import {type ChangeEvent, type SubmitEvent, useEffect, useState} from "react";
import Form from "react-bootstrap/Form";
import Button from "react-bootstrap/esm/Button";
import {apiFetch} from "../api.ts";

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
        const { name, value } = event.target;

        if (name === 'categoryId') {
            const selected = categories.find(category => String(category.id) === value);
            setRequest(prev => ({
                ...prev,
                categoryId: value === '' ? null : value,
                category: selected?.name ?? '',
            }));
            return;
        }

        setRequest(prev => ({ ...prev, [name]: value }));
    }

    return (
        <>
            <h1>Create Lot</h1>
            <Form noValidate onSubmit={handleSubmit}>
                <Form.Group className="mb-3" controlId="form-name">
                    <Form.Label>Email</Form.Label>
                    <Form.Control
                        type="name"
                        name="name"
                        onChange={handleChange}
                        value={request.name ?? ''}
                    />
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-description">
                    <Form.Label>Email</Form.Label>
                    <Form.Control
                        type="description"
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
                <Button variant="outline-secondary" type="button">Сохранить черновик</Button>{' '}
                <Button variant="primary" type="submit">Сохранить и опубликовать</Button>
            </Form>
        </>
    )
}

export default CreateLot;