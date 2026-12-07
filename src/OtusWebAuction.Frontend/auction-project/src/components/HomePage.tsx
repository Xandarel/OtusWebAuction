import {Component} from "react";
import Showcase from './Showcase.tsx'

class HomePage extends Component
{
    render() {
        return <>
            <section>
                <h1>Аукцион</h1>
                <Showcase />
            </section>
        </>
    }
}

export default HomePage;