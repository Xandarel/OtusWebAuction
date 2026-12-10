import {type ChangeEvent, type SubmitEvent, useEffect, useState} from "react";
import Form from "react-bootstrap/Form";
import Button from "react-bootstrap/esm/Button";
import {apiFetch} from "../api.ts";
import DatePicker from "react-datepicker";
import "react-datepicker/dist/react-datepicker.css";
import decimalRegex from "./validation.ts"

interface LotProps {
    name: string | null;
    description: string | null;
    category : string | null;
    categoryId: string | null;
    startPrice: number| null;
    buyoutPrice: number | null;
    minStep: number | null;
    endAt: Date | null;
}

interface LotError{
    responceError: string|null;
}

interface CategoryDto {
    id: number;
    name: string;
}

function CreateLot(){
    const  [request, setRequest] = useState<LotProps>({
        name: '',
        description: '',
        category: '',
        categoryId: null,
        startPrice: 0,
        buyoutPrice: 0,
        minStep: 0,
        endAt: null
    });
    const [categories, setCategories] = useState<CategoryDto[]>([]);
    const [categoriesError, setCategoriesError] = useState<string | null>(null);

    useEffect(() => {
        async function loadCategories() {
            try {
                const response = await apiFetch('/Category/GetAllPerentCategory');
                if (!response.ok) {
                    setCategoriesError('Не удалось загрузить категории');
                    return;
                }
                const data: CategoryDto[] = await response.json();
                setCategories(data);
            } catch {
                setCategoriesError('Сервер недоступен');
            }
        }

        void loadCategories();
    }, []);

    async function handleSubmit(event: SubmitEvent<HTMLFormElement>): Promise<void> {

    }

    function handleChange(event: ChangeEvent<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>) {
        const  name = event.target.name;
        let value = event.target.value;
        const char = value[value.length - 1]; // последний введённый символ

        if (char && !isValidChar(char)) {
            value = value.slice(0, -1);
        }

        if (name === 'categoryId') {
            const selected = categories.find(category => String(category.id) === value);
            setRequest(prev => ({
                ...prev,
                categoryId: value === '' ? null : value,
                category: selected?.name ?? '',
            }));
            return;
        }
        else if (name === 'endAt') {
            setRequest(prev => ({
                ...prev,
                endAt: value === '' ? null : new Date(value),
            }));
            return;
        }
        else if (name === 'startPrice')
        {
            setRequest(prev => ({
                ...prev,
                [name]: value === '' ? null : Number(value),
            }));
            setRequest(prev => ({
                ...prev,
                ['buyoutPrice']: value === '' ? null : Number(value),
            }));
            return;
        }
        else if (name === 'buyoutPrice' || name === 'minStep') {
            setRequest(prev => ({
                ...prev,
                [name]: value === '' ? null : Number(value),
            }));
            return;
        }
        else {
            setRequest(prev => ({ ...prev, [name]: value }));
        }
    }

    function toDateTimeLocalValue(date: Date | null): string {
        if (date === null) {
            return '';
        }

        const pad = (part: number) => String(part).padStart(2, '0');
        return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
    }

    function isValidChar(char: string): boolean {
        return decimalRegex.test(char);
    }

    return (
        <>
            <h1>Create Lot</h1>
            <Form noValidate onSubmit={handleSubmit}>
                <Form.Group className="mb-3" controlId="form-name">
                    <Form.Label>Название</Form.Label>
                    <Form.Control
                        type="text"
                        name="name"
                        onChange={handleChange}
                        value={request.name ?? ''}
                    />
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-description">
                    <Form.Label>Описание лота</Form.Label>
                    <Form.Control
                        as="textarea"
                        rows={3}
                        type="text"
                        name="description"
                        onChange={handleChange}
                        value={request.description ?? ''}
                    />
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-category">
                    <Form.Label>Категория</Form.Label>
                    <Form.Select
                        name="categoryId"
                        value={request.categoryId ?? ''}
                        onChange={handleChange}
                    >
                        <option value="">Выберите категорию</option>
                        {categories.map(category => (
                            <option key={category.id} value={category.id}>
                                {category.name}
                            </option>
                        ))}
                    </Form.Select>
                    {categoriesError !== null && <Form.Text className="text-danger">{categoriesError}</Form.Text>}
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-name">
                    <Form.Label>Стартовая цена</Form.Label>
                    <Form.Control
                        type="number"
                        min={0}
                        step="0.01"
                        name="startPrice"
                        onChange={handleChange}
                        value={request.startPrice ?? ''}
                    />
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-name">
                    <Form.Label>Цена выкупа лота</Form.Label>
                    <Form.Control
                        type="number"
                        min={0}
                        step="0.01"
                        name="buyoutPrice"
                        onChange={handleChange}
                        value={request.buyoutPrice ?? ''}
                    />
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-name">
                    <Form.Label>Минимальный шаг ставки</Form.Label>
                    <Form.Control
                        type="number"
                        min={0}
                        step="0.01"
                        name="minStep"
                        onChange={handleChange}
                        value={request.minStep ?? ''}
                    />
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-end-at">
                    <Form.Label>Окончание торгов</Form.Label>
                    <DatePicker
                        selected={request.endAt}
                        onChange={(date: Date | null) =>
                            setRequest(prev => ({ ...prev, endAt: date }))
                        }
                        showTimeSelect
                        timeFormat="HH:mm"
                        timeIntervals={15}
                        dateFormat="dd.MM.yyyy HH:mm"
                        minDate={new Date()}
                        placeholderText="Выберите дату и время"
                        className="form-control"
                        wrapperClassName="d-block w-100"
                    />
                </Form.Group>
                <Button variant="outline-secondary" name="draft" type="submit">
                    Сохранить черновик
                </Button>{' '}
                <Button variant="primary" type="submit" name="publish">
                    Сохранить и опубликовать
                </Button>
            </Form>
        </>
    )
}

export default CreateLot;